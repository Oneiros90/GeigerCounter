using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// @kurtdekker - Geiger Counter simulator
//
// To use:
//	- make a new scene with AudioListener (the one on the Camera will suffice)
// 	- drop this script on a blank GameObject
//	- make a UI.Slider
//		- if you don't then you will need to call DriveChance yourself
public class GeigerAudioTicker : MonoBehaviour
{
    public class Tick
    {
        public float Amplitude;
        public float Phase;
    }

    private readonly List<Tick> _ticks = new();

    [SerializeField, Range(0f, 1f)]
    private float _intensity;
    
    [SerializeField]
    private float _gain = 0.5F;
    
    [SerializeField]
    private AnimationCurve _powerCurve = AnimationCurve.Linear(0, 0, 1, 1);

    // radiation... it's all around you every day
    private const float BackgroundRadiation = 0.000001f;

    // and this is when you stick your head in the nuclear furnace
    private const float Span = 0.0100f;
    private const int NumStoredRandoms = 256000;

    private bool _running;
    private float _chance;
    private int _randomRover;
    private float[] _storedRandoms;
    private float _outputSampleRate;

    public float Intensity
    {
        get => _intensity;
        set => _intensity = value;
    }

    private IEnumerator Start()
    {
        _chance = BackgroundRadiation;

        _storedRandoms = new float[NumStoredRandoms];
        for (var i = 0; i < NumStoredRandoms; i++)
        {
            _storedRandoms[i] = Random.value;
        }

        gameObject.AddComponent<AudioSource>();

        _running = true;

        // refresh the random source to keep it new and exciting for the ear
        var fillRover = 0;
        while (true)
        {
            _outputSampleRate = AudioSettings.outputSampleRate;
            
            for (var i = 0; i < NumStoredRandoms / 50; i++)
            {
                _storedRandoms[fillRover] = Random.value;
                fillRover++;
                if (fillRover >= _storedRandoms.Length)
                {
                    fillRover = 0;
                }
            }

            yield return null;
        }
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (!_running)
        {
            return;
        }

        var dataLen = data.Length / channels;
        
        var power = _powerCurve.Evaluate(_intensity);
        power *= 44100f / _outputSampleRate;
        _chance = BackgroundRadiation + Span * power;

        var n = 0;
        while (n < dataLen)
        {
            // render all the ongoing ticks
            foreach (var tick in _ticks)
            {
                var x = _gain * tick.Amplitude * Mathf.Sin(tick.Phase);
                var i = 0;

                // random extra idea: might be kinda fun to have each
                // tick also track its left / right stereo position,
                // so that the ticks seem to come from everywhere...
                //
                // Volume wise:
                // To do this you'd need to choose and store $channels
                // worth of overall gain levels per tick and use them
                // here when writing the samples into a stream.
                //
                // Phase error wise:
                // I think if each Tick stored a phase error and used
                // it to render a second x sample above for left/right

                while (i < channels)
                {
                    data[n * channels + i] += x;
                    i++;
                }

                tick.Phase += tick.Amplitude * 0.3f;
                tick.Amplitude *= 0.993f;
            }

            // did an ionizing radiation event occur this sample frame?
            var v = _storedRandoms[_randomRover];
            if (v < _chance)
            {
                var tick = new Tick
                {
                    Amplitude = 1.0f
                };
                _ticks.Add(tick);
            }

            _randomRover++;
            if (_randomRover >= _storedRandoms.Length)
            {
                _randomRover = 0;
            }

            n++;
        }

        // tidy up lazily when ticks get pretty quiet
        _ticks.RemoveAll(x => x.Amplitude < 0.01f);
    }
}